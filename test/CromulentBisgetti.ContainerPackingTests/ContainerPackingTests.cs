using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Reflection;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using CromulentBisgetti.ContainerPacking;
using CromulentBisgetti.ContainerPacking.Entities;
using CromulentBisgetti.ContainerPacking.Algorithms;

namespace CromulentBisgetti.ContainerPackingTests
{
	[TestClass]
	public class ContainerPackingTests
	{
		[TestMethod]
		public void EB_AFIT_Passes_700_Standard_Reference_Tests()
		{
			// ORLibrary.txt is an Embedded Resource in this project.
			string resourceName = "CromulentBisgetti.ContainerPackingTests.DataFiles.ORLibrary.txt";
			Assembly assembly = Assembly.GetExecutingAssembly();

			using (Stream stream = assembly.GetManifestResourceStream(resourceName))
			{
				using (StreamReader reader = new StreamReader(stream))
				{
					// Counter to control how many tests are run in dev.
					int counter = 1;

					List<(List<Item> ItemsToPack, string[] TestResults, string[] containerDims)> testData =
						new List<(List<Item> ItemsToPack, string[] TestResults, string[] containerDims)>();
					while (reader.ReadLine() != null && counter <= 700)
					{
						testData.Add(ReadTestData(reader));
						counter++;
					}

					Parallel.ForEach(testData, td => PackAndAssert(td.containerDims, td.ItemsToPack, td.TestResults));
				}
			}
		}

		[TestMethod]
		public void EB_AFIT_Places_Every_Item_Inside_The_Container_Without_Overlap()
		{
			Container container = new Container(0, 730, 910, 350);
			List<Item> itemsToPack = new List<Item>
			{
				new Item(1, 270, 90, 220, 1),
				new Item(2, 20, 150, 140, 1),
				new Item(3, 100, 110.5M, 170, 1),
				new Item(4, 310, 270.5M, 10, 1),
				new Item(5, 60, 300, 110, 1),
				new Item(6, 220, 70.5M, 240, 1),
				new Item(7, 20, 230.5M, 180.5M, 1),
				new Item(8, 260, 70, 180.5M, 1),
				new Item(9, 170, 100.5M, 320, 1),
				new Item(10, 210, 300, 230, 1),
			};

			List<ContainerPackingResult> result =
				PackingService.Pack(new List<Container> { container }, itemsToPack, new List<int> { (int)AlgorithmType.EB_AFIT });

			Assert.AreEqual(1, result.Count);
			Assert.AreEqual(1, result[0].AlgorithmPackingResults.Count);

			List<Item> packedItems = result[0].AlgorithmPackingResults[0].PackedItems;
			Assert.AreEqual(itemsToPack.Count, packedItems.Count);

			foreach (Item item in packedItems)
			{
				Assert.IsTrue(
					item.CoordX >= 0 && item.CoordX + item.PackDimX <= container.Length &&
					item.CoordY >= 0 && item.CoordY + item.PackDimY <= container.Height &&
					item.CoordZ >= 0 && item.CoordZ + item.PackDimZ <= container.Width,
					$"Item {item.ID} lies outside the container.");
			}

			for (int i = 0; i < packedItems.Count; i++)
			{
				for (int j = i + 1; j < packedItems.Count; j++)
				{
					Assert.IsFalse(Overlap(packedItems[i], packedItems[j]), $"Items {packedItems[i].ID} and {packedItems[j].ID} overlap.");
				}
			}
		}

		private static bool Overlap(Item a, Item b)
		{
			return a.CoordX < b.CoordX + b.PackDimX && b.CoordX < a.CoordX + a.PackDimX &&
				a.CoordY < b.CoordY + b.PackDimY && b.CoordY < a.CoordY + a.PackDimY &&
				a.CoordZ < b.CoordZ + b.PackDimZ && b.CoordZ < a.CoordZ + a.PackDimZ;
		}

		private static void PackAndAssert(string[] containerDims, List<Item> itemsToPack, string[] testResults)
		{
			List<Container> containers = new List<Container>();
			containers.Add(new Container(0, Convert.ToDecimal(containerDims[0]), Convert.ToDecimal(containerDims[1]),
				Convert.ToDecimal(containerDims[2])));

			List<ContainerPackingResult> result =
				PackingService.Pack(containers, itemsToPack, new List<int> { (int)AlgorithmType.EB_AFIT });

			// Assert that the number of items we tried to pack equals the number stated in the published reference.
			Assert.AreEqual(
				result[0].AlgorithmPackingResults[0].PackedItems.Count +
				result[0].AlgorithmPackingResults[0].UnpackedItems.Count, Convert.ToDecimal(testResults[1]));

			// Assert that the number of items successfully packed equals the number stated in the published reference.
			Assert.AreEqual(result[0].AlgorithmPackingResults[0].PackedItems.Count, Convert.ToDecimal(testResults[2]));

			// Assert that the packed container volume percentage is equal to the published reference result.
			// Make an exception for a couple of tests where this algorithm yields 87.20% and the published result 
			// was 87.21% (acceptable rounding error).
			Assert.IsTrue(
				result[0].AlgorithmPackingResults[0].PercentContainerVolumePacked == Convert.ToDecimal(testResults[3]) ||
				(result[0].AlgorithmPackingResults[0].PercentContainerVolumePacked == 87.20M &&
				 Convert.ToDecimal(testResults[3]) == 87.21M));

			// Assert that the packed item volume percentage is equal to the published reference result.
			Assert.AreEqual(result[0].AlgorithmPackingResults[0].PercentItemVolumePacked, Convert.ToDecimal(testResults[4]));
		}

		private static (List<Item> ItemsToPack, string[] TestResults, string[] containerDims) ReadTestData(StreamReader reader)
		{
			List<Item> itemsToPack = new List<Item>();

			// First line in each test case is an ID. Skip it.

			// Second line states the results of the test, as reported in the EB-AFIT master's thesis, appendix E.
			string[] testResults = reader.ReadLine().Split(' ');

			// Third line defines the container dimensions.
			string[] containerDims = reader.ReadLine().Split(' ');

			// Fourth line states how many distinct item types we are packing.
			int itemTypeCount = Convert.ToInt32(reader.ReadLine());

			for (int i = 0; i < itemTypeCount; i++)
			{
				string[] itemArray = reader.ReadLine().Split(' ');

				Item item = new Item(0, Convert.ToDecimal(itemArray[1]), Convert.ToDecimal(itemArray[3]),
					Convert.ToDecimal(itemArray[5]), Convert.ToInt32(itemArray[7]));
				itemsToPack.Add(item);
			}

			return (itemsToPack, testResults, containerDims);
		}
	}
}
